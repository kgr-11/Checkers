using Checkers;
using Microsoft.VisualBasic.Devices;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Checkers.GA
{
    public class Computer
    {
        Network computer;
        public bool IsReady;//будет готов, когда обучится
        public Computer()
        {
            IsReady = false;
            computer = new Network(new List<int> { 32, 40, 10, 1 });
        }

        //функция запуска ГА
        public void LearningNetwork()
        {
            List<int> scelet = new List<int> { 32, 40, 10, 1 };//получили размер этой сети
            //обучаем сеть генетическим алгоритмом
            int countIndivid = 15;//кол-во особей в поколении
            int countGeneration = 30;//кол-во поколений
            computer = Genetic_Algorithm.GA(scelet, countIndivid, countGeneration);
            IsReady = true;
        }

        public bool NextStepComputer(Service service,out string step_text)
        {
            // 1. получаем все возможные ходы
            var possibleStep = service.All_Possible_Move();//шашки, которыми сейчас можно сходить
            if (possibleStep.Count == 0)
            {
                step_text = "";
                return true;
            }
            // 2. выбираем лучший ход из возможных
            //key - пара: key- индекс шашки которой можно сходить, value - индекс хода из массива ходов этой шашкой
            //value - оценка этого хода
            Dictionary<KeyValuePair<Node, int>, KeyValuePair<double, int>> Scores
                = new Dictionary<KeyValuePair<Node, int>, KeyValuePair<double, int>>();//оценки каждого хода из possibleStep
                                                                                       //перебор возможных ходов
                                                                                      //здесь кроме оценки запоминаем еще, насколько шашек текущего игрока стало меньше, если он сделает такой ход
                                                                                       // т.е. пытаемся оценить, съедят нас или нет
            foreach (var Checker in possibleStep)
            {
                for (int j = 0; j < Checker.Value.Count; j++)
                {
                    var path = Checker.Value[j];
                    /*//создаем копию доски - изменяя ее, никак не изменим исходную доску
                    var copy_game_place = Service.CopyGamePlace(service.game_place);*/
                    var copy = copy_board(service.game_place);
                    int countBlack = service.CountBlack;
                    int countWhite = service.CountWhite;
                    CurrentStep currentStep = service.current_step;
                    //делаем ход на исходной доске
                    Service.MakeMove(service.game_place, path, service.current_step);
                    //преобразуем доску в список 
                    var cond = Genetic_Algorithm.Condition(service.game_place);
                    //делаем прямой проход
                    var sc = computer.Forward(cond);//получаем оценку этого хода

                    //здесь должен быть перебор ходов соперника
                    //у него надо будет выбрать лучший ход
                    // и потом запомнить, сколько шашек осталось 
                    service.ChangePace();//смена хода на ход соперника
                    StepOpponent(service);
                    //смотрим сколько осталось наших шашек - шашек текущего игрока
                    int diff=service.current_step==CurrentStep.White?countWhite-service.CountWhite:countBlack-service.CountBlack;
                    Scores[new KeyValuePair<Node, int>(Checker.Key, j)] = new KeyValuePair<double, int>(sc,diff);//запоминаем оценку
                    //откат доски до изначальной
                    service.BackLastCondition(copy, countWhite, countBlack, currentStep);
                }
            }
            //находим лучший ход
            var bestMove = Scores
                .OrderBy(pair => pair.Value.Value)   // сначала по value.value по возрастания кол-во съеденных
                .ThenByDescending(pair => pair.Value.Key)      // при равенстве — по value.key тоже по убыванию оценки
                .Select(pair => pair.Key)                      // берём ключ: (Node, int) — какой шашкой и какой ход
                .FirstOrDefault();

            // 3. делаем ход
            //делаем окончательный ход на игровой доске
            var IsWasKill = service.MakeMove(possibleStep[bestMove.Key][bestMove.Value],out step_text);
            service.ResetPossibleStep();
            //если был килл - надо проверить, вдруг еще можно срубить
            if (IsWasKill)
            {
                //запоминаем, куда поставлена шашка
                int indexFin = possibleStep[bestMove.Key][bestMove.Value].Count - 1;
                Node finishPos = possibleStep[bestMove.Key][bestMove.Value][indexFin];
                if (service.IsFinishStep(finishPos))//если больше доступных киллов нет, то смена 
                {
                    //смена хода
                    // 4. конце смена хода
                    service.ChangePace();
                    return true;
                }
                return false;
            }
            else//если килла не было, то сразу смена
            {
                //смена хода
                // 4. конце смена хода
                service.ChangePace();
                return true;
            }
        }

        int[,] copy_board(Node[,] game_place)
        {
            int[,] copy = new int[game_place.GetLength(0),game_place.GetLength(1)];
            for (int i = 0; i < copy.GetLength(0); i++)
            {
                for (int j = 0; j < copy.GetLength(1); j++)
                {
                    copy[i, j] = game_place[i, j].Value;
                }
            }
            return copy;
        }
        void StepOpponent(Service service)
        {
            bool flag = true;
            while (flag)
            {
                // 1. получаем все возможные ходы
                var possibleStep = service.All_Possible_Move();//шашки, которыми сейчас можно сходить
                if (possibleStep.Count == 0)
                    return;
                // 2. выбираем лучший ход из возможных
                //key - пара: key- индекс шашки которой можно сходить, value - индекс хода из массива ходов этой шашкой
                //value - оценка этого хода
                Dictionary<KeyValuePair<Node, int>, double> Scores
                    = new Dictionary<KeyValuePair<Node, int>, double>();//оценки каждого хода из possibleStep
                                                                        //перебор возможных ходов
                                                                        //здесь кроме оценки запоминаем еще, насколько шашек текущего игрока стало меньше, если он сделает такой ход
                                                                        // т.е. пытаемся оценить, съедят нас или нет
                foreach (var Checker in possibleStep)
                {
                    for (int j = 0; j < Checker.Value.Count; j++)
                    {
                        var path = Checker.Value[j];
                        //создаем копию доски - изменяя ее, никак не изменим исходную доску
                        var copy_game_place = Service.CopyGamePlace(service.game_place);
               
                        //делаем ход на исходной доске
                        Service.MakeMove(copy_game_place, path, service.current_step);
                        //преобразуем доску в список 
                        var cond = Genetic_Algorithm.Condition(service.game_place);
                        //делаем прямой проход
                        var sc = computer.Forward(cond);//получаем оценку этого хода
                 
                        Scores[new KeyValuePair<Node, int>(Checker.Key, j)] = sc;//запоминаем оценку
                    }
                }
                //находим лучший ход
                var minKey = Scores
                             .OrderBy(pair => pair.Value)      // Сортируем по значению
                             .Select(pair => pair.Key)         // Берем только ключи
                             .FirstOrDefault();                // Берем первый (самый минимальный)
                                                               //на этом этапе знаем пару индексов = какой шашкой ходить и какой именно ход ей делать

                // 3. делаем ход
                //делаем окончательный ход на игровой доске
                var IsWasKill = service.MakeMove(possibleStep[minKey.Key][minKey.Value],out string text);
                service.ResetPossibleStep();
                //если был килл - надо проверить, вдруг еще можно срубить
                if (IsWasKill)
                {
                    //запоминаем, куда поставлена шашка
                    int indexFin = possibleStep[minKey.Key][minKey.Value].Count - 1;
                    Node finishPos = possibleStep[minKey.Key][minKey.Value][indexFin];
                    if (service.IsFinishStep(finishPos))//если больше доступных киллов нет, то смена 
                    {
                        //смена хода
                        // 4. конце смена хода
                        service.ChangePace();
                        flag = false;
                    }
                }
                else//если килла не было, то сразу смена
                {
                    //смена хода
                    // 4. конце смена хода
                    service.ChangePace();
                    flag = false;
                }
            }
        }
    }

}