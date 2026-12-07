using Microsoft.VisualBasic.Devices;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Checkers.GA
{
    public static class Genetic_Algorithm
    {
        public static Network GA(List<int> scelet, int countIndivid, int countGeneration)
        {
            Random random = new Random();

            //генерация начальной популяции
            List<KeyValuePair<Network, int>> Population = new List<KeyValuePair<Network, int>>();
            for (int i = 0; i < countIndivid; i++)
            {
                Population.Add(new KeyValuePair<Network, int>(new Network(scelet), 0));//генерация особей популяции c нулевым рейтингом
            }

            //контейнер для элитных особей
            List<KeyValuePair<Network, int>> elites = new List<KeyValuePair<Network, int>>();
            
            //идем по поколениям
            for (int generation = 0; generation <= countGeneration; generation++)
            {
                Console.WriteLine($"Поколение: {generation+1}");
                // каждое поколение к популяции добавляются 15 новых сетей
                for (int _ = 0; _ < 15; _++)
                {
                    Population.Add(new KeyValuePair<Network, int>(new Network(scelet), 0));
                }
                //Console.WriteLine("Начало турнирного отбора");
                //турнирный отбор - селекция
                for(int i=0;i<Population.Count;i++)
                {
                    //Console.WriteLine($"Играет сеть: {i + 1}");
                    Network net = Population[i].Key;
                    //сеть играет 5 игр подряд со случайными противниками одним цветом
                    HashSet<Network> opponents=new HashSet<Network>();
                    for (int _ = 0; _ < 5; _++)
                    { 
                        int index_opp=random.Next(0, Population.Count);
                        if (opponents.Contains(Population[index_opp].Key) || Population[index_opp].Key == net)
                        {
                            _--;
                            continue;
                        }
                        Network opponent = Population[index_opp].Key;
                        //игра
                        var result = Competition(net,opponent);
                        if (result == net)  //  победила первая сеть
                        {
                            Population[i] = new KeyValuePair<Network, int>(net, Population[i].Value + 1);
                            Population[index_opp] = new KeyValuePair<Network, int>(opponent, Population[index_opp].Value - 2);
                        }
                        else if (result == opponent)  // победила вторая сеть
                        {
                            Population[i] = new KeyValuePair<Network, int>(net, Population[i].Value -2);
                            Population[index_opp] = new KeyValuePair<Network, int>(opponent, Population[index_opp].Value +1);
                        }

                        //запоминаем с кем играли
                        opponents.Add(opponent);
                    }
                }
                //Console.WriteLine("Конец турнирного отбора");
                //применение элитизма
                //Console.WriteLine("Начало элитизма");
                //  сортируем популяцию по рейтингу и 15 особей с наибольшим рейтингом добавляем в контейнер
                elites = Population.OrderByDescending(x => x.Value).Take(15).ToList();
                if (generation == countGeneration)
                    break;
                //Console.WriteLine("Конец элитизма");
                //Console.WriteLine("Начало скрещивания");
                //скрещивание
                // создаем особей после мутации - сейчас сохраняем их в виде набора хромосом
                List<List<double>> newPopulation = new List<List<double>>();
                double chance = 1; //скрещиваются все между собой, никто не проталкивается дальше, только элита
                for (int k = 0; k < Population.Count(); k += 2)
                {
                    //два рандомных родителя, т.к. селекция была рандомной
                    int index1 = k;
                    int index2 = k + 1;
                    //их наборы хромосом
                    var coll1 = Population[index1].Key.chromosomes;
                    var coll2 = Population[index2].Key.chromosomes;
                    if (random.NextDouble() > chance)//клонирование двух родителей
                    {
                        newPopulation.Add(new List<double>(coll1));
                        newPopulation.Add(new List<double>(coll2));
                        continue;
                    }
                    //скрещивание 
                    List<double> newColl1 = new List<double>();
                    List<double> newColl2 = new List<double>();
                    //идем по генам - выбираем кому из потомков отдать ген первого предка, кому второго
                    for (int i = 0; i < coll1.Count(); i++)
                    {
                        if (random.Next(0, 2) == 0)
                        {
                            newColl1.Add(coll1[i]);
                            newColl2.Add(coll2[i]);
                        }
                        else
                        {
                            newColl1.Add(coll2[i]);
                            newColl2.Add(coll1[i]);
                        }
                    }
                    //формируем потомков
                    newPopulation.Add(newColl1);
                    newPopulation.Add(newColl2);
                }
                //Console.WriteLine("Конец скрещивания");
                //Console.WriteLine("Начало мутации");
                //мутации
                double persectageMutations = 0.30;//30% особей мутируют
                chance = 0.1;//10% генов мутируют
                for (int k = 0; k < newPopulation.Count(); k++)
                {
                    if (random.NextDouble() > persectageMutations)//особь не мутирует
                        continue;
                    //если мутирует, то изменяем ее гены, ! но не все, а какой-то процент
                    for (int j = 0; j < newPopulation[k].Count(); j++)
                    {
                        if (random.NextDouble() < chance)//ген мутируем
                        {
                            if (random.Next(0, 2) == 1)//+0.5
                            {
                                newPopulation[k][j] += 0.5;
                            }
                            else//-0.5
                            {
                                newPopulation[k][j] -= 0.5;
                            }
                        }
                    }
                }
                //Console.WriteLine("Конец мутации");
                //сохранение новой популяции
                Population.Clear();//очищаем текущую популяцию
                //Замена популяции на countIndivid - 15 потомков и 15 элитных
                HashSet<int>indexInPopulation= new HashSet<int>();  
                for (int _ = 0; _ < countIndivid - elites.Count(); _++)
                {
                    int index = random.Next(0, newPopulation.Count);
                    if (indexInPopulation.Contains(index))
                    {
                        _--;
                        continue;
                    }
                    Population.Add(new KeyValuePair<Network, int>(new Network(scelet, newPopulation[index]), 0));
                    indexInPopulation.Add(index);
                }
                //рандомно в популяцию вставляем элитных особей
                for (int i = 0; i < elites.Count(); i++)
                {
                    int indexInsert = random.Next(0, Population.Count());
                    Population.Insert(indexInsert, new KeyValuePair<Network, int>(elites[i].Key, 0));
                }
                Console.WriteLine($"Рейтинг самой элитной: {elites.OrderByDescending(x => x.Value).Take(1).ToList()[0].Value}");
                Console.WriteLine($"Конец поколения: {generation+1}");
            }
            //возвращаем самую элитную особь
            return Population.OrderByDescending(x => x.Value).Take(1).ToList()[0].Key;
        }

        private static Network? Competition(Network WhiteNet, Network BlackNet)
        {
            //создаем сервис игры
            Service service = new Service();

            var currNetwork = WhiteNet;
            //сети начинают играть
            int count = 0;
            while (true)
            {
                // 1. получаем все возможные ходы
                var possibleStep = service.All_Possible_Move();//шашки, которыми сейчас можно сходить
                if (possibleStep.Count == 0)//победил соперник
                {
                    if (currNetwork == WhiteNet)//сейчас ходят белые, а ходов нет - победили черные
                    {
                        return BlackNet;
                    }
                    else  //сейчас ходят черные, а ходов нет -> победили белые
                    {
                        return WhiteNet;
                    }
                }
               /* if (currNetwork == WhiteNet)
                    Console.WriteLine($"Ход белых, осталось, белых: {service.CountWhite}, черных: {service.CountBlack}");
                else
                    Console.WriteLine($"Ход черных, осталось, белых: {service.CountWhite}, черных: {service.CountBlack}");*/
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
                        var sc = currNetwork.Forward(cond);//получаем оценку этого хода

                        //здесь должен быть перебор ходов соперника
                        //у него надо будет выбрать лучший ход
                        // и потом запомнить, сколько шашек осталось 
                        service.ChangePace();//смена хода на ход соперника
                        //перебираем ходы соперника
                        StepOpponent(service,currNetwork==WhiteNet?BlackNet:WhiteNet);
                        //смотрим сколько осталось наших шашек - шашек текущего игрока
                        int diff = service.current_step == CurrentStep.White ? countWhite - service.CountWhite : countBlack - service.CountBlack;
                        Scores[new KeyValuePair<Node, int>(Checker.Key, j)] = new KeyValuePair<double, int>(sc, diff);//запоминаем оценку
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
                var IsWasKill = service.MakeMove(possibleStep[bestMove.Key][bestMove.Value], out string text);
                service.ResetPossibleStep();
                //если был килл - надо проверить, вдруг еще можно срубить
                if (IsWasKill)
                {
                    //запоминаем, куда поставлена шашка
                    int indexFin = possibleStep[bestMove.Key][bestMove.Value].Count - 1;
                    Node finishPos = possibleStep[bestMove.Key][bestMove.Value][indexFin];
                    if (service.IsFinishStep(finishPos))//если больше доступных киллов нет, то смена 
                    {
                        // 4. конце смена хода
                        service.ChangePace();
                        currNetwork = currNetwork == WhiteNet ? BlackNet : WhiteNet;
                    }
                    count++;
                }
                else//если килла не было, то сразу смена
                {
                    // 4. конце смена хода
                    service.ChangePace();
                    currNetwork = currNetwork == WhiteNet ? BlackNet : WhiteNet;
                    count++;
                }

                if (count >= 50)// если 15 ходов без взятия -> ничья
                {
                    return null;
                }
            }
            return null;
        }
        static int[,] copy_board(Node[,] game_place)
        {
            int[,] copy = new int[game_place.GetLength(0), game_place.GetLength(1)];
            for (int i = 0; i < copy.GetLength(0); i++)
            {
                for (int j = 0; j < copy.GetLength(1); j++)
                {
                    copy[i, j] = game_place[i, j].Value;
                }
            }
            return copy;
        }
        public static List<double> Condition(Node[,] game_place)
        {
            List<double> currentCondition = new List<double>();//текущее состояние
            for (int i = 0; i < game_place.GetUpperBound(0) + 1; i++)
            {
                for (int j = 0; j < game_place.GetUpperBound(1) + 1; j++)
                {
                    if ((j + 1) % 2 == 0 && (i + 1) % 2 != 0 || (j + 1) % 2 != 0 && (i + 1) % 2 == 0)
                    {
                        currentCondition.Add(game_place[i, j].Value);
                    }
                }
            }
            return currentCondition;
        }
        static void StepOpponent(Service service,Network computer)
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
                var IsWasKill = service.MakeMove(possibleStep[minKey.Key][minKey.Value], out string text);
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